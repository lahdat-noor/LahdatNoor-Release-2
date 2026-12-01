# Lahdat Noor — Release 2

Lahdat Noor (لحظة نور) is an Arabic augmented reality (AR) assistive system developed to support Deaf and Hard-of-Hearing (DHH) worshippers during congregational prayers. It combines a Unity-based mobile application with XREAL Beam Pro and XREAL Air 2 Pro smart glasses to display verified Quranic text and visual prayer guidance based on the Imam's recitation and prayer movements.

## Key Features

- **Verified Quranic Text Display:** Tracks the Imam's recitation and displays corresponding Quranic text from a verified database, with word-level synchronization and controlled recovery mechanisms.
- **Prayer Movement Guidance:** Displays visual cues for prayer transitions, including bowing (Ruku'), prostration (Sujud), and other supported prayer states.
- **Mosque Discovery and Broadcast Access:** Allows worshippers to search for supported mosques, manage favorites, and join active broadcasts.
- **Accessibility Settings:** Supports customization of Quranic text size and color on the smart glasses.
- **Imam Prayer Management:** Supports prayer schedules, recitation plans, manual broadcasts, and automatic broadcasting for the five daily obligatory prayers.
- **Sequential Reading and Ramadan Khatmah:** Helps Imams plan Quranic readings across rak'ahs and distribute recitation across selected prayers during Ramadan.
- **Announcements and Notifications:** Supports mosque announcements, scheduled publication, and configurable prayer reminders.
- **Administration:** Allows administrators to review mosque registration requests and manage supported mosques.
- **Listening Mode:** Provides an additional mode for displaying surrounding Arabic speech on the smart glasses without joining a mosque broadcast.

## How It Works

The system captures audio directly from the Imam through an external microphone and processes it using two complementary speech recognition paths:

- **Quranic Recitation:** NVIDIA NeMo FastConformer generates recognition results. The Quran Locator and Word Cursor mechanisms identify the corresponding position in a verified Quranic database, track word-level progression, and apply controlled recovery when recognition evidence is incomplete.
- **Prayer-Related Speech:** Microsoft Azure Speech recognizes supported prayer cues and eligible speech, including progressive Qunoot supplication transcription in supported night-prayer contexts.

The backend processes the recognition results and publishes validated Quranic text, prayer movement updates, and applicable speech captions through Supabase Realtime.

The worshipper application receives and validates these updates before presenting them through the XREAL smart glasses.

## Technologies Used

- Unity and C#
- XREAL Beam Pro and XREAL Air 2 Pro
- Python and FastAPI
- NVIDIA NeMo FastConformer
- Microsoft Azure Speech
- Supabase (Authentication, Database, and Realtime)
- Firebase Cloud Messaging (FCM)

## Project Scope

The system supports Arabic and is currently focused on supported mosques in Riyadh, Saudi Arabia. Its prayer scope includes the five daily obligatory prayers, Taraweeh, and Qiyam.

Automatic broadcast initiation is currently limited to the five daily obligatory prayers. Live broadcasting and server-based speech processing require an internet connection.

## Opening the Unity Project

1. Clone this repository with Git LFS enabled.
2. Add the cloned project folder to Unity Hub.
3. Open the project using the Unity Editor version specified in [ProjectSettings/ProjectVersion.txt](ProjectSettings/ProjectVersion.txt).

The backend server is maintained in a separate repository, linked below. Running the complete system requires its backend and cloud services to be configured.

## Backend and Project Management

- [Backend Source Code — GitHub](https://github.com/lahdat-noor/Server)
- [Backend Server — Hugging Face Spaces](https://huggingface.co/spaces/lahdat-noor-team/lahdat-noor-quran-server)
- [Jira Project Backlog](https://lahdatnoor.atlassian.net/jira/software/projects/SCRUM/boards/1/backlog)
