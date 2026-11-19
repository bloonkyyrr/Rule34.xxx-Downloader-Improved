package com.jkjakub1.r34downloader.data

import java.util.Date

/** Port of the desktop DownloadLogEntry model. */
class DownloadLogEntry {
    var id: String? = null
    var type: String? = null
    var status: String? = null
    var duration: Double = 0.0
    var fileSizeMB: Double = 0.0
    var timestamp: Date = Date()

    constructor()

    constructor(id: String?, type: String?, status: String?, duration: Double, fileSizeMB: Double = 0.0) {
        this.id = id
        this.type = type
        this.status = status
        this.duration = duration
        this.fileSizeMB = fileSizeMB
        this.timestamp = Date()
    }
}

/** Port of DownloadLogService: in-memory history of this session. */
object DownloadLogService {

    private val logs = mutableListOf<DownloadLogEntry>()

    fun addLog(id: String?, type: String?, status: String?, duration: Double, fileSizeMB: Double = 0.0) {
        synchronized(logs) {
            logs.add(DownloadLogEntry(id, type, status, duration, fileSizeMB))
        }
    }

    fun getAllLogs(): List<DownloadLogEntry> = synchronized(logs) { logs.toList() }

    fun getLogCount(): Int = synchronized(logs) { logs.size }

    fun clearLogs() {
        synchronized(logs) { logs.clear() }
    }
}
